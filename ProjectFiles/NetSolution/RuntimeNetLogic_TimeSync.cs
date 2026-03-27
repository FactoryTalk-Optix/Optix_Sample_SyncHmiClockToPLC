/*

Author:         Furio  Buonopane (GoTC)
Date:           09/06/2024

Description:    this script is used to sync time between PLC and HMI.

Note:           It is better to synchronize all program times using 'SetSystemTime' because directly setting the system time can cause various errors.
                By centralizing time synchronization through a dedicated function like SetSystemTime, you can avoid these potential pitfalls 
                and maintain the reliability and stability of your program.

*/
#region Using directives
using System;
using UAManagedCore;
using FTOptix.HMIProject;
using FTOptix.NetLogic;
using FTOptix.RAEtherNetIP;
using FTOptix.CommunicationDriver;
using System.Threading.Tasks;
using System.Threading;
#endregion

public class RuntimeNetLogic_TimeSync : BaseNetLogic
{
    public override void Start()
    {
            
     myPeriodicTask = new PeriodicTask(SetTimeFromPLC, 200, LogicObject);
     myPeriodicTask.Start();

    }
    

    public override void Stop()
    {
        
     myPeriodicTask.Dispose();
        
    }
    
    public void SetTimeFromPLC() //get PLC time and write into HMI System time
    {

        // Get variables from PLC, set the path in UI using the propertis of the script
        var present = Project.Current.GetVariable("CommDrivers/RAEtherNet_IPDriver1/RAEtherNet_IPStation1/StationStatusVariables/Synchronized");
        if ((bool)present.Value == true)

        {
            try
            {
                if (LogicObject.GetVariable("year").Value == 0)

                    // wait 5s only first time
                    Thread.Sleep(5000);

                var target = InformationModel.GetVariable(LogicObject.GetVariable("DateTimePLC").Value);
                target.RemoteRead(1000);


                int year = (Int32)LogicObject.GetVariable("year").Value;
                int month = (Int32)LogicObject.GetVariable("month").Value;
                int day = (Int32)LogicObject.GetVariable("day").Value;
                int hour = (Int32)LogicObject.GetVariable("hour").Value;
                int minute = (Int32)LogicObject.GetVariable("minute").Value;
                int second = (Int32)LogicObject.GetVariable("second").Value;

                Log.Info(year.ToString() + " " + month.ToString() + " " + day.ToString() + " " + hour.ToString() + " " + minute.ToString() + " " + second.ToString());

                // Set new time in HMI, all program that need time are link to this variable ("SetSystemTime") 
                LogicObject.GetVariable("SetHMITime").Value = new DateTime(year, month, day, hour, minute, second);
            }
            catch (Exception e)
            {

                Log.Info(e.Message);
            }
            
}
      

    }

    [ExportMethod] // Use to expose function and make it avaible from HMI UI
    public void SetTimeToPLC() // Take a variable from HMI and write into PLC to set time
    {
        // Get the variable from HMI and send to PLC
        DateTime date = LogicObject.GetVariable("SetPLCTime").Value;

        LogicObject.GetVariable("SetYear").Value = date.Year;
        LogicObject.GetVariable("SetMonth").Value = date.Month;
        LogicObject.GetVariable("SetDay").Value = date.Day;
        LogicObject.GetVariable("SetHour").Value = date.Hour;
        LogicObject.GetVariable("SetMinute").Value = date.Minute;
        LogicObject.GetVariable("SetSecond").Value = 0.0; // IT WORK'S. No need to set seconds, but without it there is a problem in the array lenght, need more investigation.

        Project.Current.GetVariable("Model/SetDateTimeCMD").Value = true; // Use the 'SetDateTimeCMD' command to change the time with a handshake. This command is designed to manage the handshake variable more effectively.

    }

    private PeriodicTask myPeriodicTask;
    private DelayedTask myDelayedTask;
}
